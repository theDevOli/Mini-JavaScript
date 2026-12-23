namespace MiniLinguagem.Compiler.Lexing;

public sealed record Token(TokenType Type, string Lexeme, int Line, int Column)
{
    /// <summary>Coluna logo após o token; é onde se aponta um ';' que faltou.</summary>
    public int EndColumn { get; init; } = Column;

    public override string ToString()
        => $"{Type,-14} '{Lexeme}' ({Line}:{Column})";
}
