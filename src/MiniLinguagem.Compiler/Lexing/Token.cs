namespace MiniLinguagem.Compiler.Lexing;

public sealed record Token(TokenType Type, string Lexeme, int Line, int Column)
{
    public override string ToString()
        => $"{Type,-14} '{Lexeme}' ({Line}:{Column})";
}
