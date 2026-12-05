using Ast.Statements;

using Lexer;

namespace Ast;

public sealed class ProgramNode : AstNode
{
    public ProgramNode(string name, BlockStatement body, SourcePosition position)
        : base(position)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(body);

        Name = name;
        Body = body;
    }

    public string Name { get; }

    public BlockStatement Body { get; }

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}