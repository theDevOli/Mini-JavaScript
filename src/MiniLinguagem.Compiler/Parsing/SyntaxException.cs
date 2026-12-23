namespace MiniLinguagem.Compiler.Parsing;

/// <summary>
/// Interrompe o comando atual do Parser. Um erro fatal interrompe a análise inteira.
/// </summary>
internal sealed class SyntaxException(string message, int line, int column, bool isFatal = false)
    : Exception(message)
{
    public int Line { get; } = line;
    public int Column { get; } = column;
    public bool IsFatal { get; } = isFatal;
}
