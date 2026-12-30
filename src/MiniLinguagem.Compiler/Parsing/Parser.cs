using MiniLinguagem.Compiler.Ast;
using MiniLinguagem.Compiler.Diagnostics;
using MiniLinguagem.Compiler.Lexing;

namespace MiniLinguagem.Compiler.Parsing;

/// <summary>
/// Analisador sintático descendente recursivo: cada produção da gramática
/// (docs/gramatica.md) corresponde a um método. Ao encontrar um erro, registra a
/// mensagem e se ressincroniza no próximo comando para continuar a análise.
/// </summary>
public sealed class Parser
{
    // Limites que impedem estouro de pilha com entradas absurdamente aninhadas.
    private const int MaxNesting = 200;
    private const int MaxOperatorsPerExpression = 1000;

    private readonly IReadOnlyList<Token> _tokens;
    private readonly DiagnosticBag _diagnostics;
    private int _current;
    private int _nesting;
    private int _operatorCount;

    public Parser(IReadOnlyList<Token> tokens, DiagnosticBag diagnostics)
    {
        _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
        _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
    }

    // programa = { comando } ;
    public ProgramNode Parse()
    {
        var statements = new List<Statement>();

        try
        {
            while (!Check(TokenType.EndOfFile))
            {
                if (Check(TokenType.RightBrace))
                {
                    ReportAt(Advance(), "'}' sem '{' correspondente.");
                    continue;
                }

                AddStatement(statements);
            }
        }
        catch (SyntaxException ex)
        {
            Report(ex);
        }

        return new ProgramNode(statements);
    }

    private void AddStatement(List<Statement> statements)
    {
        int start = _current;
        int nesting = _nesting;

        try
        {
            if (ParseStatement() is { } statement)
                statements.Add(statement);
        }
        catch (SyntaxException ex) when (!ex.IsFatal)
        {
            Report(ex);
            _nesting = nesting;
            Synchronize(start);
        }
    }

    // ----- Comandos -----

    /// <summary>Devolve <c>null</c> quando o trecho era inválido e já foi descartado.</summary>
    private Statement? ParseStatement()
    {
        switch (Peek().Type)
        {
            case TokenType.Seja:
            case TokenType.Variavel:
            case TokenType.Constante:
                return ParseDeclaration();
            case TokenType.Leia:
                return ParseRead();
            case TokenType.Escreva:
                return ParseWrite();
            case TokenType.Se:
                return ParseIf();
            case TokenType.Enquanto:
                return ParseWhile();
            case TokenType.LeftBrace:
                return ParseBlock();
            case TokenType.Identifier:
                return ParseAssignment();
            case TokenType.Senao:
                ReportAt(Advance(), "'senao' sem um 'se' correspondente.");
                return null;
            case TokenType.Semicolon:
                ReportAt(Advance(), "';' sobrando: não há comando antes dele.");
                return null;
            default:
                throw ErrorAt(Peek(), $"Esperado um comando, mas foi encontrado {Describe(Peek())}.");
        }
    }

    private DeclarationStatement? ParseDeclaration()
    {
        Token keyword = Advance();
        Token name = ExpectName($"Esperado o nome da variável depois de '{keyword.Lexeme}'");
        Expression? initializer = null;

        if (Match(TokenType.Equal))
            initializer = ParseExpression();
        else if (keyword.Type == TokenType.Constante)
        {
            ReportAt(name, $"A constante '{name.Lexeme}' precisa receber um valor na declaração.");
            // Se a linha acabou, o próximo token já é outro comando e não pode ser descartado.
            if (Peek().Line == name.Line)
                Synchronize(_current - 1);
            return null;
        }

        ExpectClosing(TokenType.Semicolon, "Faltou ';' no fim da declaração.");
        return new DeclarationStatement(keyword, name, initializer);
    }

    private AssignmentStatement? ParseAssignment()
    {
        Token name = Advance();

        if (Check(TokenType.LeftParen) || Check(TokenType.Identifier))
        {
            ReportAt(name, $"'{name.Lexeme}' não é um comando da linguagem.");
            SkipUnknownCommand();
            return null;
        }

        Expect(TokenType.Equal, $"Esperado '=' depois de '{name.Lexeme}'");
        Expression value = ParseExpression();
        ExpectClosing(TokenType.Semicolon, "Faltou ';' no fim da atribuição.");
        return new AssignmentStatement(name, value);
    }

    private ReadStatement ParseRead()
    {
        Advance();
        Expect(TokenType.LeftParen, "Esperado '(' depois de 'leia'");
        Token name = ExpectName("Esperado o nome de uma variável em 'leia'");
        ExpectClosing(TokenType.RightParen, "Faltou ')' para fechar 'leia'.");
        ExpectClosing(TokenType.Semicolon, "Faltou ';' depois de 'leia(...)'.");
        return new ReadStatement(name);
    }

    private WriteStatement ParseWrite()
    {
        Advance();
        Expect(TokenType.LeftParen, "Esperado '(' depois de 'escreva'");
        var arguments = new List<Expression>();

        if (!Check(TokenType.RightParen))
        {
            do
                arguments.Add(ParseExpression());
            while (Match(TokenType.Comma));
        }

        ExpectClosing(TokenType.RightParen, "Faltou ')' para fechar 'escreva'.");
        ExpectClosing(TokenType.Semicolon, "Faltou ';' depois de 'escreva(...)'.");
        return new WriteStatement(arguments);
    }

    private IfStatement ParseIf()
    {
        Token keyword = Advance();
        EnterNesting(keyword);

        Expression condition = ParseCondition("se");
        BlockStatement thenBranch = ParseBody("se");
        Statement? elseBranch = null;

        if (Match(TokenType.Senao))
            elseBranch = Check(TokenType.Se) ? ParseIf() : ParseBody("senao");

        _nesting--;
        return new IfStatement(condition, thenBranch, elseBranch);
    }

    private WhileStatement ParseWhile()
    {
        Advance();
        Expression condition = ParseCondition("enquanto");
        return new WhileStatement(condition, ParseBody("enquanto"));
    }

    /// <summary>
    /// Um erro dentro da condição não descarta o bloco: a análise continua a partir do '{'.
    /// </summary>
    private Expression ParseCondition(string command)
    {
        Token start = Peek();
        int nesting = _nesting;

        try
        {
            Expect(TokenType.LeftParen, $"Esperado '(' depois de '{command}'");
            Expression condition = ParseExpression();
            if (Check(TokenType.Equal))
                throw ErrorAt(Peek(), "'=' atribui um valor. Para comparar, use '=='.");
            ExpectClosing(TokenType.RightParen, $"Faltou ')' para fechar a condição de '{command}'.");
            return condition;
        }
        catch (SyntaxException ex) when (!ex.IsFatal)
        {
            Report(ex);
            _nesting = nesting;
            while (!Check(TokenType.Semicolon) && !Check(TokenType.RightBrace) && !IsAtStatementStart())
                Advance();
            return new BooleanLiteral(start);
        }
    }

    private BlockStatement ParseBody(string command)
    {
        if (Check(TokenType.LeftBrace))
            return ParseBlock();

        string message = $"Esperado '{{' depois de '{command}'";
        if (!IsAtStatementStart() && !Check(TokenType.Identifier))
            throw ErrorAt(Peek(), $"{message}, mas foi encontrado {Describe(Peek())}.");

        // Sem chaves, o comando seguinte é tratado como corpo para não gerar erros em cascata.
        ReportAfterPrevious($"{message}: o corpo precisa estar entre chaves.");
        var statements = new List<Statement>();
        EnterNesting(Peek());
        AddStatement(statements);
        _nesting--;
        return new BlockStatement(statements);
    }

    // bloco = "{", { comando }, "}" ;
    private BlockStatement ParseBlock()
    {
        Token open = Advance();
        EnterNesting(open);
        var statements = new List<Statement>();

        while (!Check(TokenType.RightBrace) && !Check(TokenType.EndOfFile))
            AddStatement(statements);

        if (!Match(TokenType.RightBrace))
            ReportAfterPrevious($"Faltou '}}' para fechar o bloco aberto na linha {open.Line}.");

        _nesting--;
        return new BlockStatement(statements);
    }

    // ----- Expressões, da menor para a maior precedência -----

    private Expression ParseExpression()
    {
        _operatorCount = 0;
        return ParseOr();
    }

    private Expression ParseOr() => ParseBinary(ParseAnd, TokenType.Ou);

    private Expression ParseAnd() => ParseBinary(ParseEquality, TokenType.E);

    private Expression ParseEquality()
        => ParseBinary(ParseRelational, TokenType.EqualEqual, TokenType.BangEqual);

    private Expression ParseRelational()
        => ParseBinary(ParseAdditive, TokenType.Greater, TokenType.Less,
            TokenType.GreaterEqual, TokenType.LessEqual);

    private Expression ParseAdditive()
        => ParseBinary(ParseMultiplicative, TokenType.Plus, TokenType.Minus);

    private Expression ParseMultiplicative()
        => ParseBinary(ParseUnary, TokenType.Star, TokenType.Slash);

    /// <summary>Produção "operando { operador operando }", associativa à esquerda.</summary>
    private Expression ParseBinary(Func<Expression> parseOperand, params TokenType[] operators)
    {
        Expression left = parseOperand();

        while (operators.Contains(Peek().Type))
        {
            Token op = Advance();
            if (++_operatorCount > MaxOperatorsPerExpression)
                throw FatalAt(op, $"Expressão grande demais: o limite é {MaxOperatorsPerExpression} operadores.");

            left = new BinaryExpression(left, op, parseOperand());
        }

        return left;
    }

    private Expression ParseUnary()
    {
        if (!Check(TokenType.Nao) && !Check(TokenType.Minus) && !Check(TokenType.Plus))
            return ParsePrimary();

        Token op = Advance();
        EnterNesting(op);
        Expression operand = ParseUnary();
        _nesting--;
        return new UnaryExpression(op, operand);
    }

    private Expression ParsePrimary()
    {
        switch (Peek().Type)
        {
            case TokenType.Number:
                return new NumberLiteral(Advance());
            case TokenType.String:
                return new StringLiteral(Advance());
            case TokenType.Verdadeiro:
            case TokenType.Falso:
                return new BooleanLiteral(Advance());
            case TokenType.Identifier:
                return new VariableExpression(Advance());
            case TokenType.LeftParen:
                EnterNesting(Advance());
                Expression expression = ParseOr();
                ExpectClosing(TokenType.RightParen, "Faltou ')' para fechar a expressão entre parênteses.");
                _nesting--;
                return expression;
            default:
                // Se a linha acabou, o erro está no fim dela, não no comando seguinte.
                if (Peek().Line > Previous().Line)
                    throw new SyntaxException($"Esperada uma expressão depois de '{Previous().Lexeme}'.",
                        Previous().Line, Previous().EndColumn);
                throw ErrorAt(Peek(), $"Esperada uma expressão, mas foi encontrado {Describe(Peek())}.");
        }
    }

    // ----- Consumo de tokens -----

    private Token Expect(TokenType type, string message)
        => Check(type)
            ? Advance()
            : throw ErrorAt(Peek(), $"{message}, mas foi encontrado {Describe(Peek())}.");

    /// <summary>
    /// Exige um nome de variável. Uma palavra reservada no lugar dele é informada e
    /// aceita como nome, para que a análise do comando continue.
    /// </summary>
    private Token ExpectName(string message)
    {
        if (!IsReservedWord(Peek().Type)
            || PeekNext().Type is not (TokenType.Equal or TokenType.Semicolon or TokenType.RightParen))
            return Expect(TokenType.Identifier, message);

        ReportAt(Peek(), $"'{Peek().Lexeme}' é uma palavra reservada e não pode ser usada como nome.");
        return Advance();
    }

    /// <summary>
    /// Exige um símbolo de fechamento (';' ou ')'). Se ele claramente só foi esquecido,
    /// registra o erro e continua como se estivesse lá.
    /// </summary>
    private void ExpectClosing(TokenType type, string message)
    {
        if (Match(type))
            return;

        bool wasForgotten = Peek().Line > Previous().Line
            || Check(TokenType.EndOfFile)
            || Check(TokenType.Semicolon)
            || Check(TokenType.RightBrace)
            || IsAtStatementStart();

        if (!wasForgotten)
            throw ErrorAt(Peek(), $"{message} Foi encontrado {Describe(Peek())}.");

        ReportAfterPrevious(message);
    }

    private bool IsAtStatementStart()
        => Peek().Type is TokenType.Seja or TokenType.Variavel or TokenType.Constante
            or TokenType.Se or TokenType.Enquanto or TokenType.Leia or TokenType.Escreva
            or TokenType.LeftBrace or TokenType.EndOfFile;

    private static bool IsReservedWord(TokenType type)
        => type is TokenType.Seja or TokenType.Variavel or TokenType.Constante
            or TokenType.Se or TokenType.Senao or TokenType.Enquanto
            or TokenType.Leia or TokenType.Escreva
            or TokenType.Verdadeiro or TokenType.Falso
            or TokenType.E or TokenType.Ou or TokenType.Nao;

    private bool Match(TokenType type)
    {
        if (!Check(type))
            return false;

        Advance();
        return true;
    }

    private bool Check(TokenType type) => Peek().Type == type;

    private Token Advance()
    {
        Token token = Peek();
        if (token.Type != TokenType.EndOfFile)
            _current++;
        return token;
    }

    private Token Peek() => _tokens[_current];

    private Token PeekNext() => _tokens[Math.Min(_current + 1, _tokens.Count - 1)];

    private Token Previous() => _tokens[Math.Max(0, _current - 1)];

    // ----- Erros e recuperação -----

    /// <summary>Avança até o provável início do próximo comando, sempre consumindo algo.</summary>
    private void Synchronize(int start)
    {
        if (_current == start)
            Advance();

        while (!IsAtStatementStart() && !Check(TokenType.RightBrace))
        {
            if (Advance().Type == TokenType.Semicolon)
                return;
        }
    }

    /// <summary>Descarta algo como <c>for (...)</c>, <c>if (...)</c> ou <c>let x = 1;</c>.</summary>
    private void SkipUnknownCommand()
    {
        int depth = 0;

        while (!Check(TokenType.EndOfFile) && !Check(TokenType.LeftBrace) && !Check(TokenType.RightBrace))
        {
            if (depth == 0 && IsAtStatementStart())
                return;

            TokenType type = Advance().Type;
            if (type == TokenType.LeftParen)
                depth++;
            else if (type == TokenType.RightParen)
                depth--;
            else if (type == TokenType.Semicolon && depth <= 0)
                return;
        }
    }

    private void EnterNesting(Token token)
    {
        if (++_nesting > MaxNesting)
            throw FatalAt(token, $"Código aninhado demais: o limite é {MaxNesting} níveis.");
    }

    private static string Describe(Token token) => token.Type switch
    {
        TokenType.EndOfFile => "o fim do arquivo",
        TokenType.String => $"o texto {TextFormatter.Quote(token.Lexeme)}",
        TokenType.Number => $"o número '{token.Lexeme}'",
        _ => $"'{token.Lexeme}'"
    };

    private static SyntaxException ErrorAt(Token token, string message)
        => new(message, token.Line, token.Column);

    private static SyntaxException FatalAt(Token token, string message)
        => new(message, token.Line, token.Column, isFatal: true);

    private void Report(SyntaxException error) => Report(error.Message, error.Line, error.Column);

    private void ReportAt(Token token, string message) => Report(message, token.Line, token.Column);

    private void ReportAfterPrevious(string message)
        => Report(message, Previous().Line, Previous().EndColumn);

    private void Report(string message, int line, int column)
    {
        // O caractere inválido já foi informado; o erro sintático da mesma linha seria só eco.
        if (!_diagnostics.HasLexicalErrorOnLine(line))
            _diagnostics.Report(DiagnosticKind.Syntactic, message, line, column);
    }
}
