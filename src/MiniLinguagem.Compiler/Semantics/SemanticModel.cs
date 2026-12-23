using MiniLinguagem.Compiler.Lexing;

namespace MiniLinguagem.Compiler.Semantics;

/// <summary>
/// Resultado da análise semântica: os símbolos e a qual deles cada nome do código se refere.
/// </summary>
public sealed class SemanticModel(IReadOnlyList<Symbol> symbols, IReadOnlyDictionary<Token, Symbol> references)
{
    public IReadOnlyList<Symbol> Symbols { get; } = symbols;

    /// <summary>O token inclui linha e coluna, portanto identifica uma única ocorrência.</summary>
    public Symbol SymbolOf(Token name) => references[name];
}
