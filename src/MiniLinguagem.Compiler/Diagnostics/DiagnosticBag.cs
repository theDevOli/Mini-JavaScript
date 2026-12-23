namespace MiniLinguagem.Compiler.Diagnostics;

/// <summary>
/// Acumula as mensagens de todas as etapas, para que uma única compilação
/// mostre todos os erros em vez de parar no primeiro.
/// </summary>
public sealed class DiagnosticBag
{
    private readonly List<Diagnostic> _items = [];

    public bool HasErrors => _items.Any(d => d.IsError);

    public void Report(DiagnosticKind kind, string message, int line, int column)
        => _items.Add(new Diagnostic(kind, message, line, column));

    public bool HasLexicalErrorOnLine(int line)
        => _items.Any(d => d.Kind == DiagnosticKind.Lexical && d.Line == line);

    public IReadOnlyList<Diagnostic> InSourceOrder()
        => _items.OrderBy(d => d.Line).ThenBy(d => d.Column).ToList();
}
