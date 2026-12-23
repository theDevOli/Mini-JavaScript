namespace MiniLinguagem.Compiler.Ast;

public static class TextFormatter
{
    /// <summary>Volta um texto já decodificado para a forma escrita no código-fonte.</summary>
    public static string Quote(string text)
        => '"' + text
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\t", "\\t") + '"';
}
