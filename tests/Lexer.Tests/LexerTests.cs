namespace Lexer.Tests;

public class LexerTests
{
    public static TheoryData<string, int, int> InvalidCharacterCases()
    {
        return new TheoryData<string, int, int>
        {
            { "a ! b", 1, 2 },
            { "a \0 b", 1, 2 },
            { "a ÿ b", 1, 2 },
            { "a\r\n?", 2, 0 },
            { "a } b", 1, 2 },
        };
    }

    [Theory]
    [MemberData(nameof(InvalidCharacterCases))]
    public void NextToken_InvalidCharacter_Throws(string sourceText, int expectedLine, int expectedColumn)
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens(sourceText));

        Assert.Equal(new SourcePosition(expectedLine, expectedColumn), ex.Position);
    }

    public static TheoryData<string, string> IdentifierCases()
    {
        return new TheoryData<string, string>
        {
            { "a", "a" },
            { "a1", "a1" },
            { "a_b", "a_b" },
            { "_a", "_a" },
            { "ABC", "abc" },
            { "begin1", "begin1" },
            { "writelnx", "writelnx" },
            { "for123", "for123" },
            { "tot", "tot" },
        };
    }

    [Theory]
    [MemberData(nameof(IdentifierCases))]
    public void NextToken_Identifier_ReturnsLowercased(string identifierText, string expectedValue)
    {
        List<Token> tokens = ScanTokens(identifierText);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal(expectedValue, tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    public static TheoryData<string, int, int> InvalidIdentifierCases()
    {
        return new TheoryData<string, int, int> { { "1a", 1, 0 }, { "абв", 1, 0 }, };
    }

    [Theory]
    [MemberData(nameof(InvalidIdentifierCases))]
    public void NextToken_InvalidIdentifier_Throws(string sourceText, int expectedLine, int expectedColumn)
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens(sourceText));

        Assert.Equal(new SourcePosition(expectedLine, expectedColumn), ex.Position);
    }

    public static TheoryData<string, TokenType> KeywordCases()
    {
        return new TheoryData<string, TokenType>
        {
            { "program", TokenType.Program },
            { "var", TokenType.Var },
            { "const", TokenType.Const },
            { "procedure", TokenType.Procedure },
            { "function", TokenType.Function },
            { "integer", TokenType.Integer },
            { "real", TokenType.Real },
            { "boolean", TokenType.Boolean },
            { "string", TokenType.String },
            { "record", TokenType.Record },
            { "array", TokenType.Array },
            { "of", TokenType.Of },
            { "begin", TokenType.Begin },
            { "end", TokenType.End },
            { "if", TokenType.If },
            { "then", TokenType.Then },
            { "else", TokenType.Else },
            { "while", TokenType.While },
            { "do", TokenType.Do },
            { "write", TokenType.Write },
            { "writeln", TokenType.Writeln },
            { "read", TokenType.Read },
            { "readln", TokenType.Readln },
            { "readreal", TokenType.ReadReal },
            { "readlnreal", TokenType.ReadlnReal },
            { "true", TokenType.True },
            { "false", TokenType.False },
            { "and", TokenType.And },
            { "or", TokenType.Or },
            { "not", TokenType.Not },
            { "div", TokenType.Div },
            { "mod", TokenType.Mod },
            { "for", TokenType.For },
            { "to", TokenType.To },
            { "break", TokenType.Break },
            { "continue", TokenType.Continue },
        };
    }

    [Theory]
    [MemberData(nameof(KeywordCases))]
    public void NextToken_Keyword_ReturnsKeyword(string keywordText, TokenType expectedType)
    {
        List<Token> tokens = ScanTokens(keywordText);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(expectedType, tokens[0].Type);
        Assert.Equal(keywordText, tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    public static TheoryData<string, TokenType> MixedCaseKeywordCases()
    {
        return new TheoryData<string, TokenType>
        {
            { "PROGRAM", TokenType.Program },
            { "Begin", TokenType.Begin },
            { "WriteLn", TokenType.Writeln },
            { "TRUE", TokenType.True },
            { "False", TokenType.False },
        };
    }

    [Theory]
    [MemberData(nameof(MixedCaseKeywordCases))]
    public void NextToken_MixedCaseKeyword_ReturnsLowercased(string keywordText, TokenType expectedType)
    {
        List<Token> tokens = ScanTokens(keywordText);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(expectedType, tokens[0].Type);
        Assert.Equal(keywordText.ToLowerInvariant(), tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    public static TheoryData<string> IntegerCases()
    {
        return
        [
            "0",
            "123",
            "2147483648",
        ];
    }

    [Theory]
    [MemberData(nameof(IntegerCases))]
    public void NextToken_Integer_ReturnsSameText(string numberText)
    {
        List<Token> tokens = ScanTokens(numberText);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.IntegerLiteral, tokens[0].Type);
        Assert.Equal(numberText, tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    public static TheoryData<string, TokenType[]> SignAndDotCases()
    {
        return new TheoryData<string, TokenType[]>
        {
            { "-1", [TokenType.Minus, TokenType.IntegerLiteral, TokenType.Eof] },
            { "-1.2", [TokenType.Minus, TokenType.RealLiteral, TokenType.Eof] },
            { "1.", [TokenType.IntegerLiteral, TokenType.Dot, TokenType.Eof] },
            { "1..5", [TokenType.IntegerLiteral, TokenType.DoubleDot, TokenType.IntegerLiteral, TokenType.Eof] },
            { "1.2/3.0", [TokenType.RealLiteral, TokenType.Slash, TokenType.RealLiteral, TokenType.Eof] },
        };
    }

    [Theory]
    [MemberData(nameof(SignAndDotCases))]
    public void NextToken_NumberWithOperators_UsesLongestTokens(string sourceText, TokenType[] expectedTokenTypes)
    {
        AssertTokenTypes(sourceText, expectedTokenTypes);
    }

    public static TheoryData<string> InvalidNumberCases() =>
    [
        "01",
        "007.5",
        "1.5e2",
        "1_"
    ];

    [Theory]
    [MemberData(nameof(InvalidNumberCases))]
    public void NextToken_InvalidNumber_Throws(string sourceText)
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens(sourceText));

        Assert.Equal(new SourcePosition(1, 0), ex.Position);
    }

    public static TheoryData<string, string> StringCases()
    {
        return new TheoryData<string, string>
        {
            { "''", string.Empty },
            { "'abc'", "abc" },
            { "'aBc'", "aBc" },
            { "'a\tb'", "a\tb" },
            { "'{}'", "{}" },
            { "'//'", "//" },
            { "'ÿ'", "ÿ" },
            { "'абв'", "абв" },
            { "'a''b'", "a'b" },
            { "''''", "'" },
        };
    }

    [Theory]
    [MemberData(nameof(StringCases))]
    public void NextToken_String_ReturnsWithoutQuotes(string sourceText, string expectedValue)
    {
        List<Token> tokens = ScanTokens(sourceText);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.StringLiteral, tokens[0].Type);
        Assert.Equal(expectedValue, tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    public static TheoryData<int> ControlCharCases()
    {
        return
        [
            0x00,
            0x0C,
            0x7F,
        ];
    }

    [Theory]
    [MemberData(nameof(ControlCharCases))]
    public void NextToken_ControlCharInString_Throws(int code)
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens("'a" + (char)code + "b'"));

        Assert.Equal(new SourcePosition(1, 2), ex.Position);
    }

    public static TheoryData<string> NextTokenUnclosedStringCases() =>
    [
        "'a\nb'", "'a\rb'", "'a", "'a''"
    ];

    [Theory]
    [MemberData(nameof(NextTokenUnclosedStringCases))]
    public void NextToken_UnclosedString_Throws(string sourceText)
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens(sourceText));

        Assert.Equal(new SourcePosition(1, 0), ex.Position);
    }

    public static TheoryData<string, TokenType> OperatorCases()
    {
        return new TheoryData<string, TokenType>
        {
            { "+", TokenType.Plus },
            { "-", TokenType.Minus },
            { "*", TokenType.Multiply },
            { "=", TokenType.Equal },
            { "<>", TokenType.NotEqual },
            { "<", TokenType.Less },
            { "<=", TokenType.LessOrEqual },
            { ">", TokenType.Greater },
            { ">=", TokenType.GreaterOrEqual },
            { ":=", TokenType.Assign },
        };
    }

    [Theory]
    [MemberData(nameof(OperatorCases))]
    public void NextToken_Operator_ReturnsOperator(string operatorText, TokenType expectedType)
    {
        List<Token> tokens = ScanTokens(operatorText);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(expectedType, tokens[0].Type);
        Assert.Equal(operatorText, tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    public static TheoryData<string, TokenType[]> AdjacentOperatorCases()
    {
        return new TheoryData<string, TokenType[]>
        {
            { ":==", [TokenType.Assign, TokenType.Equal, TokenType.Eof] },
            { "<>=", [TokenType.NotEqual, TokenType.Equal, TokenType.Eof] },
            { ": =", [TokenType.Colon, TokenType.Equal, TokenType.Eof] },
        };
    }

    [Theory]
    [MemberData(nameof(AdjacentOperatorCases))]
    public void NextToken_AdjacentOperators_UseLongestMatch(string sourceText, TokenType[] expectedTokenTypes)
    {
        AssertTokenTypes(sourceText, expectedTokenTypes);
    }

    public static TheoryData<string, TokenType> SeparatorCases()
    {
        return new TheoryData<string, TokenType>
        {
            { "(", TokenType.OpenParen },
            { ")", TokenType.CloseParen },
            { "[", TokenType.OpenBracket },
            { "]", TokenType.CloseBracket },
            { ",", TokenType.Comma },
            { ":", TokenType.Colon },
            { ";", TokenType.Semicolon },
            { ".", TokenType.Dot },
            { "..", TokenType.DoubleDot },
        };
    }

    [Theory]
    [MemberData(nameof(SeparatorCases))]
    public void NextToken_Separator_ReturnsSeparator(string separatorText, TokenType expectedType)
    {
        List<Token> tokens = ScanTokens(separatorText);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(expectedType, tokens[0].Type);
        Assert.Equal(separatorText, tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    public static TheoryData<string, TokenType[]> CodeFragmentCases()
    {
        return new TheoryData<string, TokenType[]>
        {
            { "...", [TokenType.DoubleDot, TokenType.Dot, TokenType.Eof] },
            {
                "(*a*)", [
                    TokenType.OpenParen, TokenType.Multiply, TokenType.Identifier, TokenType.Multiply,
                    TokenType.CloseParen, TokenType.Eof
                ]
            },
            {
                "a:array[1..10]of integer;", [
                    TokenType.Identifier, TokenType.Colon, TokenType.Array, TokenType.OpenBracket,
                    TokenType.IntegerLiteral, TokenType.DoubleDot, TokenType.IntegerLiteral, TokenType.CloseBracket,
                    TokenType.Of, TokenType.Integer, TokenType.Semicolon, TokenType.Eof,
                ]
            },
            {
                "const a = 1;", [
                    TokenType.Const, TokenType.Identifier, TokenType.Equal, TokenType.IntegerLiteral,
                    TokenType.Semicolon, TokenType.Eof
                ]
            },
            {
                "writeln('a');", [
                    TokenType.Writeln, TokenType.OpenParen, TokenType.StringLiteral, TokenType.CloseParen,
                    TokenType.Semicolon, TokenType.Eof
                ]
            },
        };
    }

    [Theory]
    [MemberData(nameof(CodeFragmentCases))]
    public void NextToken_CodeFragment_ReturnsTokens(string sourceText, TokenType[] expectedTokenTypes)
    {
        AssertTokenTypes(sourceText, expectedTokenTypes);
    }

    public static TheoryData<string, TokenType[]> CommentCases()
    {
        return new TheoryData<string, TokenType[]>
        {
            { "//abc", [TokenType.Eof] },
            { "//abc\na", [TokenType.Identifier, TokenType.Eof] },
            { "//abc\ra", [TokenType.Identifier, TokenType.Eof] },
            { "{\tabc\r\n}a", [TokenType.Identifier, TokenType.Eof] },
            { "{a{b}c", [TokenType.Identifier, TokenType.Eof] },
            { "//'{}абв\na", [TokenType.Identifier, TokenType.Eof] },
            { "{'//абв}a", [TokenType.Identifier, TokenType.Eof] },
            { "a{}b", [TokenType.Identifier, TokenType.Identifier, TokenType.Eof] },
        };
    }

    [Theory]
    [MemberData(nameof(CommentCases))]
    public void NextToken_Comment_IsSkipped(string sourceText, TokenType[] expectedTokenTypes)
    {
        AssertTokenTypes(sourceText, expectedTokenTypes);
    }

    [Fact]
    public void NextToken_NestedBlockComment_Throws()
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens("{a{b}c}"));

        Assert.Equal(new SourcePosition(1, 6), ex.Position);
    }

    [Fact]
    public void NextToken_UnclosedBlockComment_Throws()
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens("a\n{b"));

        Assert.Equal(2, ex.Line);
    }

    [Theory]
    [MemberData(nameof(ControlCharCases))]
    public void NextToken_ControlCharInLineComment_Throws(int code)
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens("//a" + (char)code + "b\nc"));

        Assert.Equal(new SourcePosition(1, 3), ex.Position);
    }

    [Theory]
    [MemberData(nameof(ControlCharCases))]
    public void NextToken_ControlCharInBlockComment_Throws(int code)
    {
        LexerException ex = Assert.Throws<LexerException>(() => ScanTokens("{a" + (char)code + "b}c"));

        Assert.Equal(1, ex.Line);
    }

    public static TheoryData<string> NextTokenEmptySourceCases() => ["", " \t\n\r\f\r\n"];

    [Theory]
    [MemberData(nameof(NextTokenEmptySourceCases))]
    public void NextToken_EmptySource_ReturnsEof(string sourceText)
    {
        AssertTokenTypes(sourceText, [TokenType.Eof]);
    }

    public static TheoryData<string, int, int> LineBreakCases()
    {
        return new TheoryData<string, int, int>
        {
            { "a\nb", 2, 0 }, { "a\rb", 2, 0 }, { "a\r\nb", 2, 0 }, { "{\n\n}  a", 3, 3 },
        };
    }

    [Theory]
    [MemberData(nameof(LineBreakCases))]
    public void NextToken_AfterLineBreak_HasNextLine(string sourceText, int expectedLine, int expectedColumn)
    {
        List<Token> tokens = ScanTokens(sourceText);

        Assert.Equal(new SourcePosition(expectedLine, expectedColumn), tokens[^2].Position);
    }

    [Fact]
    public void NextToken_MultilineSource_ReturnsPositions()
    {
        List<Token> tokens = ScanTokens("program a;\r\n  var b: integer;\r\nbegin end.");

        (TokenType Type, int Line, int Column)[] expected =
        [
            (TokenType.Program, 1, 0),
            (TokenType.Identifier, 1, 8),
            (TokenType.Semicolon, 1, 9),
            (TokenType.Var, 2, 2),
            (TokenType.Identifier, 2, 6),
            (TokenType.Colon, 2, 7),
            (TokenType.Integer, 2, 9),
            (TokenType.Semicolon, 2, 16),
            (TokenType.Begin, 3, 0),
            (TokenType.End, 3, 6),
            (TokenType.Dot, 3, 9),
            (TokenType.Eof, 3, 10),
        ];
        Assert.Equal(expected, tokens.Select(t => (t.Type, t.Line, t.Column)).ToArray());
    }

    [Fact]
    public void NextToken_ErrorInMiddle_ReturnsTokensBefore()
    {
        Lexer lexer = CreateLexer("a b @ c");

        Token first = lexer.NextToken();
        Token second = lexer.NextToken();
        LexerException exception = Assert.Throws<LexerException>(lexer.NextToken);

        Assert.Equal("a", first.Value);
        Assert.Equal("b", second.Value);
        Assert.Equal(new SourcePosition(1, 4), exception.Position);
    }

    [Fact]
    public void NextToken_AfterEof_ReturnsEof()
    {
        Lexer lexer = CreateLexer("a");
        lexer.NextToken();

        Token first = lexer.NextToken();
        Token second = lexer.NextToken();

        Assert.Equal(TokenType.Eof, first.Type);
        Assert.Equal(TokenType.Eof, second.Type);
    }

    [Fact]
    public void NextToken_FullProgram_NoErrors()
    {
        const string sourceText = """
                                  program a;
                                  const
                                    n = 10;
                                  var
                                    b: array[1..10] of integer;
                                    c: record d: string; e: boolean; end;
                                    i: integer;

                                  function f(x: integer): integer;
                                  begin
                                    f := x * 2 div 1 mod 3;
                                  end;

                                  begin
                                    readln(i);
                                    while (i <= n) and not (i = 5) do
                                    begin
                                      b[i] := -1;
                                      i := i + 1;
                                    end;
                                    c.d := 'a''b';
                                    c.e := true or false;
                                    if i <> 0 then writeln(f(i)) else read(i);
                                    if i >= 1 then write(c.d);
                                  end.
                                  """;

        List<Token> tokens = ScanTokens(sourceText);

        Assert.Equal(TokenType.Program, tokens[0].Type);
        Assert.Equal(TokenType.End, tokens[^3].Type);
        Assert.Equal(TokenType.Dot, tokens[^2].Type);
        Assert.Equal(TokenType.Eof, tokens[^1].Type);
        Assert.Contains(tokens, t => t.Type == TokenType.Const);
        Assert.Contains(tokens, t => t.Type == TokenType.Readln);
        Assert.Contains(tokens, t => t.Type == TokenType.Writeln);
    }

    [Fact]
    public void LexerException_WithPosition_IncludesPositionInMessage()
    {
        LexerException ex = new("error", new SourcePosition(3, 7));

        Assert.Equal(3, ex.Line);
        Assert.Equal(7, ex.Column);
        Assert.StartsWith("error", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Line = 3", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Column = 7", ex.Message, StringComparison.Ordinal);
    }

    private static List<Token> ScanTokens(string source)
    {
        Lexer lexer = CreateLexer(source);
        List<Token> tokens = [];
        while (true)
        {
            Token token = lexer.NextToken();
            tokens.Add(token);
            if (token.Type == TokenType.Eof)
            {
                return tokens;
            }
        }
    }

    private static void AssertTokenTypes(string sourceText, TokenType[] expectedTokenTypes)
    {
        List<Token> tokens = ScanTokens(sourceText);

        Assert.Equal(expectedTokenTypes.Length, tokens.Count);
        for (int i = 0; i < expectedTokenTypes.Length; i++)
        {
            Assert.Equal(expectedTokenTypes[i], tokens[i].Type);
        }
    }

    private static Lexer CreateLexer(string source)
    {
        return new Lexer(source);
    }
}