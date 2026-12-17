using System.Globalization;
using System.Text;

namespace MiniLinguagem.Compiler.Lexing;

/// <summary>
/// Converte os caracteres da Mini-Linguagem em português em tokens.
/// Não executa análise sintática nem semântica.
/// </summary>
public sealed class Lexer
{
    private readonly string _source;
    private readonly List<Token> _tokens = [];
    private int _start;
    private int _current;
    private int _line = 1;
    private int _column = 1;
    private int _startLine = 1;
    private int _startColumn = 1;

    private static readonly Dictionary<string, TokenType> Keywords = new()
    {
        ["seja"] = TokenType.Seja,
        ["variavel"] = TokenType.Variavel,
        ["constante"] = TokenType.Constante,
        ["se"] = TokenType.Se,
        ["senao"] = TokenType.Senao,
        ["enquanto"] = TokenType.Enquanto,
        ["leia"] = TokenType.Leia,
        ["escreva"] = TokenType.Escreva,
        ["verdadeiro"] = TokenType.Verdadeiro,
        ["falso"] = TokenType.Falso,
        ["e"] = TokenType.E,
        ["ou"] = TokenType.Ou,
        ["nao"] = TokenType.Nao
    };

    public Lexer(string source)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public IReadOnlyList<Token> ScanTokens()
    {
        while (!IsAtEnd())
        {
            _start = _current;
            _startLine = _line;
            _startColumn = _column;
            ScanToken();
        }

        _tokens.Add(new Token(TokenType.EndOfFile, string.Empty, _line, _column));
        return _tokens;
    }

    private void ScanToken()
    {
        char c = Advance();

        switch (c)
        {
            case ' ': case '\r': case '\t': case '\n':
                return;
            case '(': Add(TokenType.LeftParen); return;
            case ')': Add(TokenType.RightParen); return;
            case '{': Add(TokenType.LeftBrace); return;
            case '}': Add(TokenType.RightBrace); return;
            case ';': Add(TokenType.Semicolon); return;
            case ',': Add(TokenType.Comma); return;
            case '+': Add(TokenType.Plus); return;
            case '-': Add(TokenType.Minus); return;
            case '*': Add(TokenType.Star); return;

            case '/':
                if (Match('/'))
                {
                    SkipLineComment();
                    return;
                }
                if (Match('*'))
                {
                    SkipBlockComment();
                    return;
                }
                Add(TokenType.Slash);
                return;

            case '!':
                if (Match('=')) Add(TokenType.BangEqual);
                else throw Error("O operador de negação da linguagem é a palavra 'nao'.");
                return;
            case '=':
                Add(Match('=') ? TokenType.EqualEqual : TokenType.Equal);
                return;
            case '>':
                Add(Match('=') ? TokenType.GreaterEqual : TokenType.Greater);
                return;
            case '<':
                Add(Match('=') ? TokenType.LessEqual : TokenType.Less);
                return;
            case '&':
                throw Error("Operador '&' não utilizado. Use a palavra 'e'.");
            case '|':
                throw Error("Operador '|' não utilizado. Use a palavra 'ou'.");
            case '"':
                ScanString();
                return;
        }

        if (IsDigit(c))
        {
            ScanNumber();
            return;
        }

        if (IsIdentifierStart(c))
        {
            ScanIdentifier();
            return;
        }

        throw Error($"Caractere não reconhecido: '{c}'.");
    }

    private void ScanIdentifier()
    {
        while (IsIdentifierPart(Peek()))
            Advance();

        string lexeme = CurrentLexeme();
        Add(Keywords.TryGetValue(lexeme, out TokenType type)
            ? type
            : TokenType.Identifier);
    }

    private void ScanNumber()
    {
        while (IsDigit(Peek()))
            Advance();

        if (Peek() == '.' && IsDigit(PeekNext()))
        {
            Advance();
            while (IsDigit(Peek()))
                Advance();
        }

        string lexeme = CurrentLexeme();
        if (!double.TryParse(lexeme, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out _))
            throw Error($"Número inválido: '{lexeme}'.");

        Add(TokenType.Number);
    }

    private void ScanString()
    {
        var decoded = new StringBuilder();

        while (!IsAtEnd() && Peek() != '"')
        {
            char c = Advance();

            if (c == '\n')
                throw Error("Quebra de linha não permitida dentro de string.");

            if (c != '\\')
            {
                decoded.Append(c);
                continue;
            }

            if (IsAtEnd())
                throw Error("Sequência de escape incompleta na string.");

            char escaped = Advance();
            switch (escaped)
            {
                case '\\': decoded.Append('\\'); break;
                case '"': decoded.Append('"'); break;
                case 'n': decoded.Append('\n'); break;
                case 't': decoded.Append('\t'); break;
                default:
                    throw Error($"Sequência de escape inválida: '\\{escaped}'.");
            }
        }

        if (IsAtEnd())
            throw Error("Texto não terminado. Esperado '\"'.");

        Advance();
        Add(TokenType.String, decoded.ToString());
    }

    private void SkipLineComment()
    {
        while (!IsAtEnd() && Peek() != '\n')
            Advance();
    }

    private void SkipBlockComment()
    {
        while (!IsAtEnd())
        {
            if (Peek() == '*' && PeekNext() == '/')
            {
                Advance();
                Advance();
                return;
            }

            Advance();
        }

        throw Error("Comentário de bloco não terminado. Esperado '*/'.");
    }

    private void Add(TokenType type, string? value = null)
        => _tokens.Add(new Token(type, value ?? CurrentLexeme(), _startLine, _startColumn));

    private char Advance()
    {
        char c = _source[_current++];
        if (c == '\n')
        {
            _line++;
            _column = 1;
        }
        else
        {
            _column++;
        }

        return c;
    }

    private bool Match(char expected)
    {
        if (IsAtEnd() || _source[_current] != expected)
            return false;

        Advance();
        return true;
    }

    private char Peek() => IsAtEnd() ? '\0' : _source[_current];

    private char PeekNext()
        => _current + 1 >= _source.Length ? '\0' : _source[_current + 1];

    private bool IsAtEnd() => _current >= _source.Length;

    private string CurrentLexeme() => _source[_start.._current];

    private static bool IsDigit(char c) => c is >= '0' and <= '9';

    private static bool IsIdentifierStart(char c)
        => c is >= 'a' and <= 'z'
            or >= 'A' and <= 'Z'
            or '_';

    private static bool IsIdentifierPart(char c)
        => IsIdentifierStart(c) || IsDigit(c);

    private LexicalException Error(string message)
        => new(message, _startLine, _startColumn);
}
