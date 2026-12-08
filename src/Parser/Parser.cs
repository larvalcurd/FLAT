using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

namespace Parsing;

public class Parser
{
    private readonly Lexer.Lexer _lexer;
    private Token _currentToken;

    public Parser(string source)
    {
        _lexer = new Lexer.Lexer(source);
        _currentToken = _lexer.NextToken();
    }

    public ProgramNode ParseProgram()
    {
        Token program = Expect(TokenType.Program);
        Token name = Expect(TokenType.Identifier);
        Expect(TokenType.Semicolon);
        List<Declaration> declarations = ParseVariableSection();
        BlockStatement body = ParseBlock();
        Expect(TokenType.Dot);
        Expect(TokenType.Eof);

        return new ProgramNode(name.Value, declarations, body, program.Position);
    }

    private List<Declaration> ParseVariableSection()
    {
        List<Declaration> declarations = [];
        if (_currentToken.Type != TokenType.Var)
        {
            return declarations;
        }

        Advance();
        do
        {
            Token name = Expect(TokenType.Identifier);
            declarations.Add(new VariableDeclaration(name.Value, name.Position));
            while (_currentToken.Type == TokenType.Comma)
            {
                Advance();
                name = Expect(TokenType.Identifier);
                declarations.Add(new VariableDeclaration(name.Value, name.Position));
            }

            Expect(TokenType.Colon);
            Expect(TokenType.Integer);
            Expect(TokenType.Semicolon);
        }
        while (_currentToken.Type == TokenType.Identifier);

        return declarations;
    }

    private BlockStatement ParseBlock()
    {
        Token begin = Expect(TokenType.Begin);
        List<Statement> statements = [];
        while (_currentToken.Type != TokenType.End && _currentToken.Type != TokenType.Eof)
        {
            statements.Add(ParseInstruction());
            Expect(TokenType.Semicolon);
        }

        Expect(TokenType.End);
        return new BlockStatement(statements, begin.Position);
    }

    private Statement ParseInstruction()
    {
        return _currentToken.Type switch
        {
            TokenType.Write => ParseWrite(TokenType.Write, false),
            TokenType.Writeln => ParseWrite(TokenType.Writeln, true),
            TokenType.Identifier => ParseAssignment(),
            _ => throw new ParserException(
                $"Expected Write, Writeln or an assignment, found {_currentToken.Type}", _currentToken.Position),
        };
    }

    private AssignmentStatement ParseAssignment()
    {
        Token name = Expect(TokenType.Identifier);
        Expect(TokenType.Assign);
        return new AssignmentStatement(name.Value, ParseExpression(), name.Position);
    }

    private WriteStatement ParseWrite(TokenType keyword, bool appendNewLine)
    {
        Token token = Expect(keyword);
        Expect(TokenType.OpenParen);
        Expression value = ParseExpression();
        Expect(TokenType.CloseParen);

        return new WriteStatement(value, appendNewLine, token.Position);
    }

    private Expression ParseExpression()
    {
        Expression left = ParseSimpleExpression();
        BinaryOperation? operation = _currentToken.Type switch
        {
            TokenType.Equal => BinaryOperation.Equal,
            TokenType.NotEqual => BinaryOperation.NotEqual,
            TokenType.Less => BinaryOperation.LessThan,
            TokenType.LessOrEqual => BinaryOperation.LessThanOrEqual,
            TokenType.Greater => BinaryOperation.GreaterThan,
            TokenType.GreaterOrEqual => BinaryOperation.GreaterThanOrEqual,
            _ => null,
        };

        if (operation is null)
        {
            return left;
        }

        Token token = Advance();
        Expression right = ParseSimpleExpression();
        return new BinaryOperationExpression(
            left,
            operation.Value,
            right,
            token.Position
        );
    }

    private Expression ParseSimpleExpression()
    {
        Expression left = ParseTerm();
        while (true)
        {
            BinaryOperation? operation = _currentToken.Type switch
            {
                TokenType.Plus => BinaryOperation.Add,
                TokenType.Minus => BinaryOperation.Subtract,
                TokenType.Or => BinaryOperation.Or,
                _ => null,
            };

            if (operation is null)
            {
                return left;
            }

            Token token = Advance();
            Expression right = ParseTerm();
            left = new BinaryOperationExpression(
                left,
                operation.Value,
                right,
                token.Position
            );
        }
    }

    private Expression ParseTerm()
    {
        Expression left = ParseFactor();
        while (true)
        {
            BinaryOperation? operation = _currentToken.Type switch
            {
                TokenType.Multiply => BinaryOperation.Multiply,
                TokenType.Div => BinaryOperation.Divide,
                TokenType.Mod => BinaryOperation.Modulo,
                TokenType.And => BinaryOperation.And,
                _ => null,
            };

            if (operation is null)
            {
                return left;
            }

            Token token = Advance();
            Expression right = ParseFactor();
            left = new BinaryOperationExpression(
                left,
                operation.Value,
                right,
                token.Position
            );
        }
    }

    private Expression ParseFactor()
    {
        UnaryOperation? operation = _currentToken.Type switch
        {
            TokenType.Minus => UnaryOperation.Negate,
            TokenType.Not => UnaryOperation.Not,
            _ => null,
        };

        if (operation is null)
        {
            return ParsePrimary();
        }

        Token token = Advance();
        Expression operand = ParseFactor();
        return new UnaryOperationExpression(
            operation.Value,
            operand,
            token.Position
        );
    }

    private Expression ParsePrimary()
    {
        switch (_currentToken.Type)
        {
            case TokenType.OpenParen:
                Expect(TokenType.OpenParen);
                Expression expression = ParseExpression();
                Expect(TokenType.CloseParen);
                return expression;
            case TokenType.Read:
                return ParseRead(TokenType.Read);
            case TokenType.Readln:
                return ParseRead(TokenType.Readln);
            case TokenType.Identifier:
                return ParseIdentifierExpression();
        }

        Token number = Expect(TokenType.IntegerLiteral);
        if (!int.TryParse(number.Value, out int value))
        {
            throw new ParserException("Integer is out of range", number.Position);
        }

        return new LiteralExpression(value, number.Position);
    }

    private FunctionCallExpression ParseRead(TokenType keyword)
    {
        Token token = Expect(keyword);
        Expect(TokenType.OpenParen);
        Expect(TokenType.CloseParen);

        return new FunctionCallExpression(token.Value, [], token.Position);
    }

    private Expression ParseIdentifierExpression()
    {
        Token name = Expect(TokenType.Identifier);
        if (_currentToken.Type != TokenType.OpenParen)
        {
            return new VariableAccessExpression(name.Value, name.Position);
        }

        Advance();
        List<Expression> arguments = ParseExpressionList();
        Expect(TokenType.CloseParen);

        return new FunctionCallExpression(name.Value, arguments, name.Position);
    }

    private List<Expression> ParseExpressionList()
    {
        List<Expression> arguments = [ParseExpression()];
        while (_currentToken.Type == TokenType.Comma)
        {
            Expect(TokenType.Comma);
            arguments.Add(ParseExpression());
        }

        return arguments;
    }

    private Token Expect(TokenType expected)
    {
        return _currentToken.Type != expected
            ? throw new ParserException($"Expected {expected}, found {_currentToken.Type}", _currentToken.Position)
            : Advance();
    }

    private Token Advance()
    {
        Token token = _currentToken;
        _currentToken = _lexer.NextToken();
        return token;
    }
}