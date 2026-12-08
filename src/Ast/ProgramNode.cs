using Ast.Declarations;
using Ast.Statements;

using Lexer;

namespace Ast;

public sealed class ProgramNode : AstNode
{
    public ProgramNode(string name, List<Declaration> declarations, BlockStatement body, SourcePosition position)
        : base(position)
    {
        Name = name;
        Declarations = declarations;
        Body = body;
    }

    public string Name { get; }

    public List<Declaration> Declarations { get; }

    public BlockStatement Body { get; }

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}