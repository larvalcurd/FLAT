using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

namespace Semantics.Passes;

public sealed class CheckTypesPass : AbstractPass
{
    public override void Visit(AssignmentStatement node)
    {
        base.Visit(node);
        CheckType(node.Value, node.Variable!.DeclaredType, "Assignment value");
    }

    public override void Visit(VariableDeclaration node)
    {
        base.Visit(node);
        if (node.DefaultValue is not null)
        {
            CheckType(node.DefaultValue, node.DeclaredType, "Default value");
        }
    }

    public override void Visit(ReturnStatement node)
    {
        base.Visit(node);
        if (node.Value is not null)
        {
            CheckType(node.Value, node.Subprogram!.ReturnType, "Return value");
        }
    }

    public override void Visit(IfElseStatement node)
    {
        base.Visit(node);
        CheckType(node.Condition, DataType.Boolean, "If condition");
    }

    public override void Visit(WhileLoopStatement node)
    {
        base.Visit(node);
        CheckType(node.Condition, DataType.Boolean, "While condition");
    }

    public override void Visit(ForLoopStatement node)
    {
        base.Visit(node);
        CheckType(node.Counter!.DeclaredType, DataType.Integer, "For counter", node.CounterPosition);
        CheckType(node.StartValue, DataType.Integer, "For start value");
        CheckType(node.EndValue, DataType.Integer, "For end value");
    }

    private static void CheckType(Expression value, DataType? expected, string subject)
    {
        CheckType(value.ResultType, expected, subject, value.Position);
    }

    private static void CheckType(DataType? actual, DataType? expected, string subject, SourcePosition position)
    {
        if (actual != expected)
        {
            throw new SemanticException($"{subject} must have type {expected}, got {actual}", position);
        }
    }
}