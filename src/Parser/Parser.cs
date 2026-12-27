using System.Runtime.CompilerServices;

using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using MicroPascal;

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
        List<Declaration> declarations = [.. ParseVariableSection()];
        while (_currentToken.Type is TokenType.Function or TokenType.Procedure)
        {
            declarations.Add(ParseFunctionDeclaration());
        }

        BlockStatement body = ParseBlock();
        Expect(TokenType.Dot);
        Expect(TokenType.Eof);

        return new ProgramNode(name.Value, declarations, body, program.Position);
    }

    private List<VariableDeclaration> ParseVariableSection()
    {
        List<VariableDeclaration> declarations = [];
        if (_currentToken.Type != TokenType.Var)
        {
            return declarations;
        }

        Advance();
        do
        {
            ParseVariableDeclarations(declarations);
            Expect(TokenType.Semicolon);
        }
        while (_currentToken.Type == TokenType.Identifier);

        return declarations;
    }

    private void ParseVariableDeclarations(List<VariableDeclaration> declarations)
    {
        List<Token> names = [Expect(TokenType.Identifier)];
        while (_currentToken.Type == TokenType.Comma)
        {
            Advance();
            names.Add(Expect(TokenType.Identifier));
        }

        Expect(TokenType.Colon);
        DataType type = ParseType();
        foreach (Token name in names)
        {
            declarations.Add(new VariableDeclaration(name.Value, name.Position, type));
        }
    }

    private DataType ParseType()
    {
        DataType type = _currentToken.Type switch
        {
            TokenType.Integer => DataType.Integer,
            TokenType.Real => DataType.Real,
            TokenType.Boolean => DataType.Boolean,
            _ => throw new ParserException(
                $"Expected Integer, Real or Boolean, found {_currentToken.Type}", _currentToken.Position),
        };
        Advance();
        return type;
    }

    private FunctionDeclaration ParseFunctionDeclaration()
    {
        Token keyword = Advance();
        Token name = Expect(TokenType.Identifier);
        List<VariableDeclaration> parameters = ParseParameterDeclarationList();
        DataType? returnType = null;
        if (keyword.Type == TokenType.Function)
        {
            Expect(TokenType.Colon);
            returnType = ParseType();
        }

        Expect(TokenType.Semicolon);
        List<VariableDeclaration> localVariables = ParseVariableSection();
        BlockStatement body = ParseBlock();
        Expect(TokenType.Semicolon);

        return new FunctionDeclaration(
            name.Value,
            returnType,
            parameters,
            localVariables,
            body,
            name.Position
        );
    }

    private List<VariableDeclaration> ParseParameterDeclarationList()
    {
        Expect(TokenType.OpenParen);
        List<VariableDeclaration> parameters = [];
        if (_currentToken.Type != TokenType.CloseParen)
        {
            ParseParameterDeclarations(parameters);
            while (_currentToken.Type == TokenType.Semicolon)
            {
                Advance();
                ParseParameterDeclarations(parameters);
            }
        }

        Expect(TokenType.CloseParen);
        return parameters;
    }

    private void ParseParameterDeclarations(List<VariableDeclaration> parameters)
    {
        List<Token> names = [Expect(TokenType.Identifier)];
        while (_currentToken.Type == TokenType.Comma)
        {
            Advance();
            names.Add(Expect(TokenType.Identifier));
        }

        Expect(TokenType.Colon);
        DataType type = ParseType();
        Expression? defaultValue = null;
        if (_currentToken.Type == TokenType.Equal)
        {
            Token equalToken = Advance();
            if (names.Count > 1)
            {
                throw new ParserException(
                    "Default value is only allowed for a single parameter",
                    equalToken.Position);
            }

            defaultValue = ParseDefaultValue();
        }

        foreach (Token name in names)
        {
            parameters.Add(new VariableDeclaration(name.Value, name.Position, type, defaultValue));
        }
    }

    private Expression ParseDefaultValue()
    {
        SourcePosition pos = _currentToken.Position;
        bool isNegative = false;

        if (_currentToken.Type == TokenType.Minus)
        {
            isNegative = true;
            Advance();
        }

        switch (_currentToken.Type)
        {
            case TokenType.True or TokenType.False:
                {
                    if (isNegative)
                    {
                        throw new ParserException("Default value cannot be negative for boolean type", pos);
                    }

                    Token boolean = Advance();
                    return new LiteralExpression(boolean.Type == TokenType.True, pos);
                }

            case TokenType.IntegerLiteral:
                {
                    Token number = Advance();
                    return !int.TryParse(number.Value, out int value) ? throw new ParserException("Integer is out of range", number.Position) : new LiteralExpression(isNegative ? -value : value, pos);
                }

            case TokenType.RealLiteral:
                {
                    Token real = Advance();
                    return !RealNumber.TryParse(real.Value, out float valueReal) ? throw new ParserException("Real is out of range", real.Position) : new LiteralExpression(isNegative ? -valueReal : valueReal, pos);
                }

            default:
                throw new ParserException(
                    $"Expected a literal as default value, found {_currentToken.Type}",
                    _currentToken.Position);
        }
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
        RuntimeHelpers.EnsureSufficientExecutionStack();
        return _currentToken.Type switch
        {
            TokenType.Begin => ParseBlock(),
            TokenType.If => ParseIf(),
            TokenType.While => ParseWhile(),
            TokenType.For => ParseFor(),
            TokenType.Break => new BreakStatement(Advance().Position),
            TokenType.Continue => new ContinueStatement(Advance().Position),
            TokenType.Write => ParseWrite(TokenType.Write, false),
            TokenType.Writeln => ParseWrite(TokenType.Writeln, true),
            TokenType.Return => ParseReturn(),
            TokenType.Identifier => ParseIdentifierStatement(),
            _ => throw new ParserException(
                $"Expected a statement, found {_currentToken.Type}", _currentToken.Position),
        };
    }

    private IfElseStatement ParseIf()
    {
        Token keyword = Expect(TokenType.If);
        Expression condition = ParseExpression();
        Expect(TokenType.Then);
        Statement thenBranch = ParseInstruction();
        Statement? elseBranch = null;
        if (_currentToken.Type == TokenType.Else)
        {
            Advance();
            elseBranch = ParseInstruction();
        }

        return new IfElseStatement(condition, thenBranch, elseBranch, keyword.Position);
    }

    private WhileLoopStatement ParseWhile()
    {
        Token keyword = Expect(TokenType.While);
        Expression condition = ParseExpression();
        Expect(TokenType.Do);
        return new WhileLoopStatement(condition, ParseInstruction(), keyword.Position);
    }

    private ForLoopStatement ParseFor()
    {
        Token keyword = Expect(TokenType.For);
        Token counter = Expect(TokenType.Identifier);
        Expect(TokenType.Assign);
        Expression start = ParseExpression();
        Expect(TokenType.To);
        Expression end = ParseExpression();
        Expect(TokenType.Do);
        return new ForLoopStatement(counter.Value, counter.Position, start, end, ParseInstruction(), keyword.Position);
    }

    private Statement ParseIdentifierStatement()
    {
        Token name = Expect(TokenType.Identifier);
        if (_currentToken.Type == TokenType.Assign)
        {
            Advance();
            return new AssignmentStatement(name.Value, ParseExpression(), name.Position);
        }

        return new CallStatement(ParseCall(name));
    }

    private ReturnStatement ParseReturn()
    {
        Token keyword = Expect(TokenType.Return);
        Expression? value = _currentToken.Type is TokenType.Semicolon or TokenType.Else ? null : ParseExpression();
        return new ReturnStatement(value, keyword.Position);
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
                TokenType.Slash => BinaryOperation.RealDivide,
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
        RuntimeHelpers.EnsureSufficientExecutionStack();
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
            case TokenType.Read or TokenType.Readln or TokenType.ReadReal or TokenType.ReadlnReal:
                return ParseRead();
            case TokenType.RealLiteral:
                Token real = Advance();
                return !RealNumber.TryParse(real.Value, out float valueReal)
                    ? throw new ParserException("Real is out of range", real.Position)
                    : new LiteralExpression(valueReal, real.Position);
            case TokenType.True or TokenType.False:
                Token boolean = Advance();
                return new LiteralExpression(boolean.Type == TokenType.True, boolean.Position);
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

    private FunctionCallExpression ParseRead()
    {
        Token token = Advance();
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

        return ParseCall(name);
    }

    private FunctionCallExpression ParseCall(Token name)
    {
        Expect(TokenType.OpenParen);
        List<Expression> arguments = _currentToken.Type == TokenType.CloseParen ? [] : ParseExpressionList();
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