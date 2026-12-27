using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

namespace Semantics.Passes;

public abstract class AbstractPass : IAstVisitor
{
    public virtual void Visit(ProgramNode node)
    {
        foreach (Declaration declaration in node.Declarations)
        {
            declaration.Accept(this);
        }

        node.Body.Accept(this);
    }

    public virtual void Visit(BlockStatement node)
    {
        foreach (Statement statement in node.Statements)
        {
            statement.Accept(this);
        }
    }

    public virtual void Visit(WriteStatement node)
    {
        node.Value.Accept(this);
    }

    public virtual void Visit(LiteralExpression node)
    {
    }

    public virtual void Visit(UnaryOperationExpression node)
    {
        node.Operand.Accept(this);
    }

    public virtual void Visit(BinaryOperationExpression node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);
    }

    public virtual void Visit(FunctionCallExpression node)
    {
        foreach (Expression argument in node.Arguments)
        {
            argument.Accept(this);
        }
    }

    public virtual void Visit(VariableDeclaration node)
    {
        node.DefaultValue?.Accept(this);
    }

    public virtual void Visit(VariableAccessExpression node)
    {
    }

    public virtual void Visit(AssignmentStatement node)
    {
        node.Value.Accept(this);
    }

    public virtual void Visit(FunctionDeclaration node)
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

    public virtual void Visit(CallStatement node)
    {
        node.Call.Accept(this);
    }

    public virtual void Visit(ReturnStatement node)
    {
        node.Value?.Accept(this);
    }

    public virtual void Visit(IfElseStatement node)
    {
        node.Condition.Accept(this);
        node.ThenBranch.Accept(this);
        node.ElseBranch?.Accept(this);
    }

    public virtual void Visit(WhileLoopStatement node)
    {
        node.Condition.Accept(this);
        VisitLoopBody(node.LoopBody);
    }

    public virtual void Visit(ForLoopStatement node)
    {
        node.StartValue.Accept(this);
        node.EndValue.Accept(this);
        VisitLoopBody(node.LoopBody);
    }

    public virtual void Visit(BreakStatement node)
    {
    }

    public virtual void Visit(ContinueStatement node)
    {
    }

    protected virtual void VisitLoopBody(Statement body)
    {
        body.Accept(this);
    }
}