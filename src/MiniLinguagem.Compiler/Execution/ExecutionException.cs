namespace MiniLinguagem.Compiler.Execution;

/// <summary>Erro que só aparece quando o programa roda, como somar um número a um texto digitado.</summary>
public sealed class ExecutionException(string message) : Exception(message);
