namespace MiniLinguagem.Compiler.Lexing;

public sealed class LexicalException : Exception
{
    public int Line { get; }
    public int Column { get; }

    public LexicalException(string message, int line, int column)
        : base($"Erro léxico na linha {line}, coluna {column}: {message}")
    {
        Line = line;
        Column = column;
    }
}
