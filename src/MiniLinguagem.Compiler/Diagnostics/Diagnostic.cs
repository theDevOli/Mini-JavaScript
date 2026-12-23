namespace MiniLinguagem.Compiler.Diagnostics;

public enum DiagnosticKind
{
    Lexical,
    Syntactic,
    Semantic,
    Warning
}

/// <summary>Mensagem do compilador ligada a uma posição do código-fonte.</summary>
public sealed record Diagnostic(DiagnosticKind Kind, string Message, int Line, int Column)
{
    public bool IsError => Kind != DiagnosticKind.Warning;

    public override string ToString()
    {
        string prefix = Kind switch
        {
            DiagnosticKind.Lexical => "Erro léxico",
            DiagnosticKind.Syntactic => "Erro sintático",
            DiagnosticKind.Semantic => "Erro semântico",
            _ => "Aviso"
        };

        return $"{prefix} na linha {Line}, coluna {Column}: {Message}";
    }
}
