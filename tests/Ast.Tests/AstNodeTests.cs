using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

namespace Ast.Tests;

public class AstNodeTests
{
    [Fact]
    public void Accept_Program_VisitsNodesInOrder()
    {
        SourcePosition position = new(1, 1);

        LiteralExpression two = new(2, position);
        UnaryOperationExpression minusTwo = new(
            UnaryOperation.Negate,
            two,
            position
        );

        FunctionCallExpression read = new(
            "read",
            [],
            new SourcePosition(3, 1)
        );
        BinaryOperationExpression sum = new(
            minusTwo,
            BinaryOperation.Add,
            read,
            position
        );
        WriteStatement write = new(
            sum,
            true,
            position
        );
        BlockStatement body = new([write], position);

        ProgramNode program = new(
            "Demo",
            [],
            body,
            position
        );
        RecordingVisitor visitor = new();

        program.Accept(visitor);

        Assert.Equal([program, body, write, sum, minusTwo, two, read], visitor.Nodes);
        Assert.Equal(new SourcePosition(3, 1), read.Position);
    }

    [Fact]
    public void Constructor_InputListsChanged_PreservesTree()
    {
        SourcePosition position = new(1, 1);

        LiteralExpression two = new(2, position);
        List<Expression> arguments = [two];

        FunctionCallExpression abs = new(
            "abs",
            arguments,
            position
        );

        WriteStatement write = new(
            abs,
            true,
            position
        );

        List<Statement> statements = [write];
        BlockStatement block = new(statements, position);

        arguments.Clear();
        statements.Clear();

        Assert.Same(two, Assert.Single(abs.Arguments));
        Assert.Same(write, Assert.Single(block.Statements));
    }

    [Fact]
    public void Clear_ReadOnlyNodeCollections_ThrowsNotSupportedException()
    {
        SourcePosition position = new(1, 1);
        FunctionCallExpression abs = new("abs", [new LiteralExpression(2, position)], position);
        BlockStatement block = new([new WriteStatement(abs, true, position)], position);

        Exception? argumentsError = Record.Exception(() => ((IList<Expression>)abs.Arguments).Clear());
        Exception? statementsError = Record.Exception(() => ((IList<Statement>)block.Statements).Clear());

        Assert.IsType<NotSupportedException>(argumentsError);
        Assert.IsType<NotSupportedException>(statementsError);
    }

    private class RecordingVisitor : IAstVisitor
    {
        public List<AstNode> Nodes { get; } = [];

        public void Visit(ProgramNode node)
        {
            Nodes.Add(node);
            foreach (Declaration declaration in node.Declarations)
            {
                declaration.Accept(this);
            }

            node.Body.Accept(this);
        }

        public void Visit(BlockStatement node)
        {
            Nodes.Add(node);
            foreach (Statement statement in node.Statements)
            {
                statement.Accept(this);
            }
        }

        public void Visit(WriteStatement node)
        {
            Nodes.Add(node);
            node.Value.Accept(this);
        }

        public void Visit(BinaryOperationExpression node)
        {
            Nodes.Add(node);
            node.Left.Accept(this);
            node.Right.Accept(this);
        }

        public void Visit(UnaryOperationExpression node)
        {
            Nodes.Add(node);
            node.Operand.Accept(this);
        }

        public void Visit(FunctionCallExpression node)
        {
            Nodes.Add(node);
            foreach (Expression argument in node.Arguments)
            {
                argument.Accept(this);
            }
        }

        public void Visit(LiteralExpression node)
        {
            Nodes.Add(node);
        }

        public void Visit(VariableDeclaration node)
        {
            Nodes.Add(node);
        }

        public void Visit(VariableAccessExpression node)
        {
            Nodes.Add(node);
        }

        public void Visit(AssignmentStatement node)
        {
            Nodes.Add(node);
            node.Value.Accept(this);
        }

        public void Visit(FunctionDeclaration node)
        {
            Nodes.Add(node);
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
            Nodes.Add(node);
            node.Call.Accept(this);
        }

        public void Visit(ReturnStatement node)
        {
            Nodes.Add(node);
            node.Value?.Accept(this);
        }

        public void Visit(IfElseStatement node)
        {
            Nodes.Add(node);
            node.Condition.Accept(this);
            node.ThenBranch.Accept(this);
            node.ElseBranch?.Accept(this);
        }

        public void Visit(WhileLoopStatement node)
        {
            Nodes.Add(node);
            node.Condition.Accept(this);
            node.LoopBody.Accept(this);
        }

        public void Visit(ForLoopStatement node)
        {
            Nodes.Add(node);
            node.StartValue.Accept(this);
            node.EndValue.Accept(this);
            node.LoopBody.Accept(this);
        }

        public void Visit(BreakStatement node)
        {
            Nodes.Add(node);
        }

        public void Visit(ContinueStatement node)
        {
            Nodes.Add(node);
        }
    }
}