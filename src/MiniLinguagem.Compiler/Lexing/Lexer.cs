using System.Globalization;
using System.Text;
using MiniLinguagem.Compiler.Diagnostics;

namespace MiniLinguagem.Compiler.Lexing;

/// <summary>
/// Converte os caracteres da Mini-Linguagem em português em tokens.
/// Não executa análise sintática nem semântica.
/// Sem <see cref="DiagnosticBag"/>, lança <see cref="LexicalException"/> no primeiro erro;
/// com ele, registra o erro, recupera-se e continua até o fim do arquivo.
/// </summary>
public sealed class Lexer
{
    private readonly string _source;
    private readonly DiagnosticBag? _diagnostics;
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

    public Lexer(string source, DiagnosticBag? diagnostics = null)
    {
        _diagnostics = diagnostics;
        _source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public IReadOnlyList<Token> ScanTokens()
    {
        while (!IsAtEnd())
        {
            _start = _current;
            _startLine = _line;
            _startColumn = _column;

            try
            {
                ScanToken();
            }
            catch (LexicalException ex) when (_diagnostics is not null)
            {
                Record(ex);
            }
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
                if (Match('='))
                {
                    Add(TokenType.BangEqual);
                    return;
                }
                Report("O operador de negação da linguagem é a palavra 'nao'.");
                Add(TokenType.Nao);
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
                Match('&');
                Report("Operador '&' não utilizado. Use a palavra 'e'.");
                Add(TokenType.E);
                return;
            case '|':
                Match('|');
                Report("Operador '|' não utilizado. Use a palavra 'ou'.");
                Add(TokenType.Ou);
                return;
            case '"':
                ScanString();
                return;
        }

        if (IsDigit(c))
        {
            ScanNumber();
            return;
        }

        if (IsIdentifierStart(c) || char.IsLetter(c))
        {
            ScanIdentifier();
            return;
        }

        throw Error($"Caractere não reconhecido: '{c}'.");
    }

    private void ScanIdentifier()
    {
        ConsumeWord();

        string lexeme = CurrentLexeme();
        if (!lexeme.All(IsIdentifierPart))
        {
            ReportAccentedWord(lexeme);
            return;
        }

        Add(Keywords.TryGetValue(lexeme, out TokenType type)
            ? type
            : TokenType.Identifier);
    }

    private void ConsumeWord()
    {
        while (IsIdentifierPart(Peek()) || char.IsLetter(Peek()))
            Advance();
    }

    /// <summary>
    /// Trata palavras como "senão": informa o erro e segue com a forma sem acento.
    /// </summary>
    private void ReportAccentedWord(string word)
    {
        string plain = RemoveAccents(word);
        bool isKeyword = Keywords.TryGetValue(plain, out TokenType type);

        Report(isKeyword
            ? $"'{word}' não é reconhecido. A palavra reservada é '{plain}', sem acento."
            : $"Identificador inválido: '{word}'. Use apenas letras sem acento, números e '_'.");
        Add(isKeyword ? type : TokenType.Identifier);
    }

    private static string RemoveAccents(string word)
        => string.Concat(word.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));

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

        if (IsIdentifierStart(Peek()) || char.IsLetter(Peek()))
        {
            ConsumeWord();
            Report($"Identificador inválido: '{CurrentLexeme()}'. Identificadores não podem começar com número.");
            Add(TokenType.Identifier);
            return;
        }

        string lexeme = CurrentLexeme();
        if (!double.TryParse(lexeme, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out double value) || double.IsInfinity(value))
            throw Error($"Número inválido: '{lexeme}'.");

        Add(TokenType.Number);
    }

    private void ScanString()
    {
        var decoded = new StringBuilder();

        while (!IsAtEnd() && Peek() != '"')
        {
            if (Peek() == '\n')
            {
                Report("Quebra de linha não permitida dentro de string. Faltou fechar as aspas?");
                Add(TokenType.String, decoded.ToString());
                return;
            }

            char c = Advance();

            if (c != '\\')
            {
                decoded.Append(c);
                continue;
            }

            if (IsAtEnd() || Peek() is '\n' or '\r')
            {
                Report("Sequência de escape incompleta na string.");
                continue;
            }

            char escaped = Advance();
            switch (escaped)
            {
                case '\\': decoded.Append('\\'); break;
                case '"': decoded.Append('"'); break;
                case 'n': decoded.Append('\n'); break;
                case 't': decoded.Append('\t'); break;
                default:
                    Report($"Sequência de escape inválida: '\\{escaped}'.");
                    break;
            }
        }

        if (IsAtEnd())
            Report("Texto não terminado. Esperado '\"'.");
        else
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
        => _tokens.Add(new Token(type, value ?? CurrentLexeme(), _startLine, _startColumn)
        {
            EndColumn = _column
        });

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

    /// <summary>Informa um erro do qual o Scanner consegue se recuperar.</summary>
    private void Report(string message)
    {
        LexicalException error = Error(message);
        if (_diagnostics is null)
            throw error;

        Record(error);
    }

    private void Record(LexicalException error)
        => _diagnostics!.Report(DiagnosticKind.Lexical, error.Detail, error.Line, error.Column);

    private LexicalException Error(string message)
        => new(message, _startLine, _startColumn);
}
